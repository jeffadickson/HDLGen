`timescale 1ns/1ps
module hdlgen_rs_demo (input wire clk, input wire rst, input wire in_valid,
    input wire [7:0] sym_in, output reg out_valid, output reg [7:0] sym_out);
    wire [7:0] prod;
    assign prod[0] = sym_in[0] ^ sym_in[5] ^ sym_in[7];
    assign prod[1] = sym_in[0] ^ sym_in[1] ^ sym_in[6];
    assign prod[2] = sym_in[1] ^ sym_in[2] ^ sym_in[5];
    assign prod[3] = sym_in[0] ^ sym_in[2] ^ sym_in[3] ^ sym_in[5] ^ sym_in[6] ^ sym_in[7];
    assign prod[4] = sym_in[1] ^ sym_in[3] ^ sym_in[4] ^ sym_in[5] ^ sym_in[6];
    assign prod[5] = sym_in[2] ^ sym_in[4] ^ sym_in[5] ^ sym_in[6] ^ sym_in[7];
    assign prod[6] = sym_in[3] ^ sym_in[5] ^ sym_in[6] ^ sym_in[7];
    assign prod[7] = sym_in[4] ^ sym_in[6] ^ sym_in[7];
    always @(posedge clk) begin if (rst) begin out_valid <= 0; sym_out <= 0; end else begin out_valid <= in_valid; sym_out <= prod; end end
endmodule
