`timescale 1ns/1ps
module hdlgen_median8_demo (input wire clk, input wire rst, input wire in_valid,
    input wire signed [15:0] in_0,
    input wire signed [15:0] in_1,
    input wire signed [15:0] in_2,
    input wire signed [15:0] in_3,
    input wire signed [15:0] in_4,
    input wire signed [15:0] in_5,
    input wire signed [15:0] in_6,
    input wire signed [15:0] in_7,
    output reg out_valid, output reg signed [15:0] median_out);
    wire signed [15:0] s0_0 = in_0;
    wire signed [15:0] s0_1 = in_1;
    wire signed [15:0] s0_2 = in_2;
    wire signed [15:0] s0_3 = in_3;
    wire signed [15:0] s0_4 = in_4;
    wire signed [15:0] s0_5 = in_5;
    wire signed [15:0] s0_6 = in_6;
    wire signed [15:0] s0_7 = in_7;
    wire signed [15:0] s1_0 = (s0_0 > s0_1) ? s0_1 : s0_0;
    wire signed [15:0] s1_1 = (s0_0 > s0_1) ? s0_0 : s0_1;
    wire signed [15:0] s1_2 = (s0_2 < s0_3) ? s0_3 : s0_2;
    wire signed [15:0] s1_3 = (s0_2 < s0_3) ? s0_2 : s0_3;
    wire signed [15:0] s1_4 = (s0_4 > s0_5) ? s0_5 : s0_4;
    wire signed [15:0] s1_5 = (s0_4 > s0_5) ? s0_4 : s0_5;
    wire signed [15:0] s1_6 = (s0_6 < s0_7) ? s0_7 : s0_6;
    wire signed [15:0] s1_7 = (s0_6 < s0_7) ? s0_6 : s0_7;
    wire signed [15:0] s2_0 = (s1_0 > s1_2) ? s1_2 : s1_0;
    wire signed [15:0] s2_2 = (s1_0 > s1_2) ? s1_0 : s1_2;
    wire signed [15:0] s2_1 = (s1_1 > s1_3) ? s1_3 : s1_1;
    wire signed [15:0] s2_3 = (s1_1 > s1_3) ? s1_1 : s1_3;
    wire signed [15:0] s2_4 = (s1_4 < s1_6) ? s1_6 : s1_4;
    wire signed [15:0] s2_6 = (s1_4 < s1_6) ? s1_4 : s1_6;
    wire signed [15:0] s2_5 = (s1_5 < s1_7) ? s1_7 : s1_5;
    wire signed [15:0] s2_7 = (s1_5 < s1_7) ? s1_5 : s1_7;
    wire signed [15:0] s3_0 = (s2_0 > s2_1) ? s2_1 : s2_0;
    wire signed [15:0] s3_1 = (s2_0 > s2_1) ? s2_0 : s2_1;
    wire signed [15:0] s3_2 = (s2_2 > s2_3) ? s2_3 : s2_2;
    wire signed [15:0] s3_3 = (s2_2 > s2_3) ? s2_2 : s2_3;
    wire signed [15:0] s3_4 = (s2_4 < s2_5) ? s2_5 : s2_4;
    wire signed [15:0] s3_5 = (s2_4 < s2_5) ? s2_4 : s2_5;
    wire signed [15:0] s3_6 = (s2_6 < s2_7) ? s2_7 : s2_6;
    wire signed [15:0] s3_7 = (s2_6 < s2_7) ? s2_6 : s2_7;
    wire signed [15:0] s4_0 = (s3_0 > s3_4) ? s3_4 : s3_0;
    wire signed [15:0] s4_4 = (s3_0 > s3_4) ? s3_0 : s3_4;
    wire signed [15:0] s4_1 = (s3_1 > s3_5) ? s3_5 : s3_1;
    wire signed [15:0] s4_5 = (s3_1 > s3_5) ? s3_1 : s3_5;
    wire signed [15:0] s4_2 = (s3_2 > s3_6) ? s3_6 : s3_2;
    wire signed [15:0] s4_6 = (s3_2 > s3_6) ? s3_2 : s3_6;
    wire signed [15:0] s4_3 = (s3_3 > s3_7) ? s3_7 : s3_3;
    wire signed [15:0] s4_7 = (s3_3 > s3_7) ? s3_3 : s3_7;
    wire signed [15:0] s5_0 = (s4_0 > s4_2) ? s4_2 : s4_0;
    wire signed [15:0] s5_2 = (s4_0 > s4_2) ? s4_0 : s4_2;
    wire signed [15:0] s5_1 = (s4_1 > s4_3) ? s4_3 : s4_1;
    wire signed [15:0] s5_3 = (s4_1 > s4_3) ? s4_1 : s4_3;
    wire signed [15:0] s5_4 = (s4_4 > s4_6) ? s4_6 : s4_4;
    wire signed [15:0] s5_6 = (s4_4 > s4_6) ? s4_4 : s4_6;
    wire signed [15:0] s5_5 = (s4_5 > s4_7) ? s4_7 : s4_5;
    wire signed [15:0] s5_7 = (s4_5 > s4_7) ? s4_5 : s4_7;
    wire signed [15:0] s6_0 = (s5_0 > s5_1) ? s5_1 : s5_0;
    wire signed [15:0] s6_1 = (s5_0 > s5_1) ? s5_0 : s5_1;
    wire signed [15:0] s6_2 = (s5_2 > s5_3) ? s5_3 : s5_2;
    wire signed [15:0] s6_3 = (s5_2 > s5_3) ? s5_2 : s5_3;
    wire signed [15:0] s6_4 = (s5_4 > s5_5) ? s5_5 : s5_4;
    wire signed [15:0] s6_5 = (s5_4 > s5_5) ? s5_4 : s5_5;
    wire signed [15:0] s6_6 = (s5_6 > s5_7) ? s5_7 : s5_6;
    wire signed [15:0] s6_7 = (s5_6 > s5_7) ? s5_6 : s5_7;
    always @(posedge clk) begin if (rst) begin out_valid <= 0; median_out <= 0; end else begin out_valid <= in_valid; median_out <= s6_4; end end
endmodule
