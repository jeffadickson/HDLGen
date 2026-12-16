`timescale 1ns/1ps
module hdlgen_crc8_demo (input wire clk, input wire rst, input wire in_valid,
    input wire [7:0] data_in, output reg [7:0] crc_out);
    wire [7:0] crc_next;
    assign crc_next[0] = crc_out[0] ^ crc_out[6] ^ crc_out[7] ^ data_in[0] ^ data_in[6] ^ data_in[7];
    assign crc_next[1] = crc_out[0] ^ crc_out[1] ^ crc_out[6] ^ data_in[0] ^ data_in[1] ^ data_in[6];
    assign crc_next[2] = crc_out[0] ^ crc_out[1] ^ crc_out[2] ^ crc_out[6] ^ data_in[0] ^ data_in[1] ^ data_in[2] ^ data_in[6];
    assign crc_next[3] = crc_out[1] ^ crc_out[2] ^ crc_out[3] ^ crc_out[7] ^ data_in[1] ^ data_in[2] ^ data_in[3] ^ data_in[7];
    assign crc_next[4] = crc_out[2] ^ crc_out[3] ^ crc_out[4] ^ data_in[2] ^ data_in[3] ^ data_in[4];
    assign crc_next[5] = crc_out[3] ^ crc_out[4] ^ crc_out[5] ^ data_in[3] ^ data_in[4] ^ data_in[5];
    assign crc_next[6] = crc_out[4] ^ crc_out[5] ^ crc_out[6] ^ data_in[4] ^ data_in[5] ^ data_in[6];
    assign crc_next[7] = crc_out[5] ^ crc_out[6] ^ crc_out[7] ^ data_in[5] ^ data_in[6] ^ data_in[7];
    always @(posedge clk) begin if (rst) crc_out <= 8'd0; else if (in_valid) crc_out <= crc_next; end
endmodule
