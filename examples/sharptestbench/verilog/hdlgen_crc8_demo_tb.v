`timescale 1ns/1ps
module hdlgen_crc8_demo_tb;
    reg clk=0, rst=1, in_valid=0; reg [7:0] data_in=0; wire [7:0] crc_out;
    always #5 clk = ~clk;
    hdlgen_crc8_demo dut(.clk(clk),.rst(rst),.in_valid(in_valid),.data_in(data_in),.crc_out(crc_out));
    initial begin
        repeat(2) @(posedge clk); rst = 0;
        @(negedge clk); in_valid = 1; data_in = 8'hA5; @(posedge clk); #1;
        if (crc_out !== 8'd114) $fatal(1);
        @(negedge clk); data_in = 8'h3C; @(posedge clk); #1;
        if (crc_out !== 8'd237) $fatal(1);
        $display("PASS: hdlgen_crc8_demo"); $finish;
    end
endmodule